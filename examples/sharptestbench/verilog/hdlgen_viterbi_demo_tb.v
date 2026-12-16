`timescale 1ns/1ps
module hdlgen_viterbi_demo_tb;
    reg clk=0, rst=1, in_valid=0, in_bit=0; wire out_valid; wire [1:0] code_out;
    always #5 clk = ~clk;
    hdlgen_viterbi_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.in_bit(in_bit),.out_valid(out_valid),.code_out(code_out));
    integer errors = 0;
    initial begin repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid=1; in_bit=1; @(posedge clk); #1; if (!out_valid || code_out !== 2'd3) errors = errors + 1;
        @(negedge clk); in_valid=1; in_bit=0; @(posedge clk); #1; if (!out_valid || code_out !== 2'd1) errors = errors + 1;
        @(negedge clk); in_valid=1; in_bit=1; @(posedge clk); #1; if (!out_valid || code_out !== 2'd0) errors = errors + 1;
        @(negedge clk); in_valid=1; in_bit=1; @(posedge clk); #1; if (!out_valid || code_out !== 2'd2) errors = errors + 1;
        @(negedge clk); in_valid=1; in_bit=0; @(posedge clk); #1; if (!out_valid || code_out !== 2'd2) errors = errors + 1;
        @(negedge clk); in_valid=1; in_bit=0; @(posedge clk); #1; if (!out_valid || code_out !== 2'd3) errors = errors + 1;
        if (errors == 0) $display("PASS: hdlgen_viterbi_demo"); else $fatal(1); $finish; end
endmodule
