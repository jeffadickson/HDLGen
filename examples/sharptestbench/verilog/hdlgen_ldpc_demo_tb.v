`timescale 1ns/1ps
module hdlgen_ldpc_demo_tb;
    reg clk = 0; reg rst = 1; reg in_valid = 0;
    reg [15:0] codeword = 0;
    wire out_valid;
    wire [7:0] syndrome;
    wire valid_codeword;
    always #5 clk = ~clk;
    hdlgen_ldpc_demo dut (.clk(clk), .rst(rst), .in_valid(in_valid), .codeword(codeword),
        .out_valid(out_valid), .syndrome(syndrome), .valid_codeword(valid_codeword));
    integer errors = 0;
    initial begin
        repeat (2) @(posedge clk); rst = 0;
        // All-zero codeword must pass parity check
        @(negedge clk); in_valid = 1; codeword = 16'd0;
        @(posedge clk); #1;
        if (!out_valid || syndrome !== 0 || !valid_codeword) begin
            $display("FAIL: zero codeword rejected syn=%b valid=%b", syndrome, valid_codeword);
            errors = errors + 1;
        end
        // Single-bit error at bit 0 must produce non-zero syndrome
        @(negedge clk); codeword = 16'd1;
        @(posedge clk); #1;
        if (!out_valid || valid_codeword) begin
            $display("FAIL: single-bit error not detected syn=%b", syndrome);
            errors = errors + 1;
        end
        if (errors == 0) $display("PASS: hdlgen_ldpc_demo (2 vectors)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule