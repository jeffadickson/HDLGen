`timescale 1ns/1ps
module hdlgen_cordic_demo_tb;
    reg clk=0, rst=1, in_valid=0;
    reg signed [15:0] x_in=0, y_in=0, z_in=0;
    wire out_valid; wire signed [15:0] x_out, y_out, z_out;
    always #5 clk = ~clk;
    hdlgen_cordic_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.x_in(x_in),.y_in(y_in),.z_in(z_in),.out_valid(out_valid),.x_out(x_out),.y_out(y_out),.z_out(z_out));
    initial begin
        repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid = 1; x_in = 1000; y_in = 0; z_in = 8192;
        @(posedge clk); @(negedge clk); in_valid = 0;
        repeat(7) @(posedge clk); #1;
        if (!out_valid || x_out !== 1172 || y_out !== 1157 || z_out !== 75) begin
            $display("FAIL: got (%0d,%0d,%0d) exp (1172,1157,75)", x_out, y_out, z_out); $fatal(1);
        end
        $display("PASS: hdlgen_cordic_demo"); $finish;
    end
endmodule