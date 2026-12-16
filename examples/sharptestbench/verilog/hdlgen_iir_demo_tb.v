`timescale 1ns/1ps
module hdlgen_iir_demo_tb;
    reg clk = 0; reg rst = 1; reg in_valid = 0;
    reg signed [15:0] x = 0;
    wire out_valid; wire signed [31:0] y;
    always #5 clk = ~clk;
    hdlgen_iir_demo dut (.clk(clk), .rst(rst), .in_valid(in_valid), .x(x), .out_valid(out_valid), .y(y));
    integer errors = 0;
    task step;
        input signed [15:0] xv;
        input signed [31:0] exp;
        begin
            @(negedge clk); in_valid = 1; x = xv;
            @(posedge clk); #1;
            if (!out_valid || y !== exp) begin
                $display("FAIL: x=%0d y=%0d expected=%0d", xv, y, exp);
                errors = errors + 1;
            end
        end
    endtask
    initial begin
        repeat (2) @(posedge clk); rst = 0;
        step(16, 64);
        step(0, 152);
        step(0, 106);
        step(0, 9);
        step(0, -18);
        step(0, -12);
        step(32, 128);
        step(-16, 243);
        step(8, 98);
        step(0, -9);
        step(0, 8);
        step(0, 3);
        if (errors == 0) $display("PASS: hdlgen_iir_demo (12 samples)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule
